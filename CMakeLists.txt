cmake_minimum_required(VERSION 3.21)
project(celestial LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_AUTOMOC ON)
set(CMAKE_AUTORCC ON)
if(NOT CMAKE_BUILD_TYPE)
  set(CMAKE_BUILD_TYPE Release)
endif()

find_package(Qt6 REQUIRED COMPONENTS Core Gui Network Qml Quick QuickControls2 DBus Test)

# Everything but main.cpp, shared by the app and the tests, so each source
# compiles once and a new file in src/ needs no line here.
file(GLOB celestial_sources CONFIGURE_DEPENDS src/*.cpp src/*.h)
list(REMOVE_ITEM celestial_sources ${CMAKE_SOURCE_DIR}/src/main.cpp)
add_library(celestial_core STATIC ${celestial_sources})
target_include_directories(celestial_core PUBLIC src)
target_link_libraries(celestial_core PUBLIC
  Qt6::Core Qt6::Gui Qt6::Network Qt6::Qml Qt6::Quick Qt6::QuickControls2 Qt6::DBus)
target_compile_options(celestial_core PUBLIC -Wall -Wextra)

add_executable(celestial src/main.cpp src/resources.qrc)
target_link_libraries(celestial PRIVATE celestial_core)

# The tests load the real Main.qml, so they carry the resources too.
enable_testing()
add_executable(celestial_tests tests/celestial_tests.cpp src/resources.qrc)
target_link_libraries(celestial_tests PRIVATE celestial_core Qt6::Test)
add_test(NAME celestial_tests COMMAND celestial_tests)
set_tests_properties(celestial_tests PROPERTIES ENVIRONMENT QT_QPA_PLATFORM=offscreen)

# `cmake --install build --prefix ~/.local` puts the app in the launcher
# before it is packaged; a package installs the same files under /usr.
include(GNUInstallDirs)
install(TARGETS celestial RUNTIME DESTINATION ${CMAKE_INSTALL_BINDIR})
install(FILES share/celestial.desktop DESTINATION ${CMAKE_INSTALL_DATADIR}/applications)
install(FILES share/celestial.svg DESTINATION ${CMAKE_INSTALL_DATADIR}/icons/hicolor/scalable/apps)
find_package(LayerShellQt REQUIRED)
target_link_libraries(celestial_core PUBLIC LayerShellQt::Interface X11 Xdamage Xfixes)
find_package(Python3 REQUIRED COMPONENTS Interpreter)
add_custom_target(pack ALL
  COMMAND ${Python3_EXECUTABLE} -m zipfile -c ${CMAKE_BINARY_DIR}/Celestial.mcpack manifest.json scripts
  WORKING_DIRECTORY ${CMAKE_SOURCE_DIR}/pack)
install(FILES ${CMAKE_BINARY_DIR}/Celestial.mcpack DESTINATION share/celestial)
add_test(NAME combos COMMAND node ${CMAKE_SOURCE_DIR}/tests/combos.mjs)
add_custom_command(OUTPUT ${CMAKE_BINARY_DIR}/cape-mod/libcelestial.so
    COMMAND bash ${CMAKE_SOURCE_DIR}/runtime/build.sh ${CMAKE_BINARY_DIR} ${CMAKE_SOURCE_DIR}/runtime
    DEPENDS runtime/cape.c runtime/build.sh)
add_custom_target(cape_mod ALL DEPENDS ${CMAKE_BINARY_DIR}/cape-mod/libcelestial.so)
add_dependencies(celestial cape_mod)
install(FILES ${CMAKE_BINARY_DIR}/cape-mod/libcelestial.so DESTINATION share/celestial/cape-mod)

find_package(LibArchive REQUIRED)
target_link_libraries(celestial_core PUBLIC LibArchive::LibArchive)
